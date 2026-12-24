"""One module per model. Each has:

VOXEL_MM  the size of one voxel in millimetres
SPACES    named boxes inside the model as (name, kind, low, high). High is not included.
          "items" is open room for belongings. "hiding" is where a case may build a secret
          compartment. The case generator does the building, the recipe only says where it fits.
build()   returns the Volume
"""
